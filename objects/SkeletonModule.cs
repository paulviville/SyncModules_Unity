#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class BoneData
{
	public string  UUID   { get; }
	public string? parent { get; }

	public BoneData ( string UUID, string? parent = null )
	{
		this.UUID   = UUID;
		this.parent = parent;
	}

	public BoneData ( Guid UUID, Guid? parent = null )
		: this( UUID.ToString( ), parent?.ToString( ) ) { }
}

public class BoneTransformData
{
	public string        UUID      { get; }
	public TransformData transform { get; }

	public BoneTransformData ( string UUID, TransformData transform )
	{
		this.UUID      = UUID;
		this.transform = transform;
	}

	public BoneTransformData ( Guid UUID, TransformData transform )
		: this( UUID.ToString( ), transform ) { }
}

/// <summary>
/// Bone hierarchy and bone transforms.
/// Legacy, kept for compatibility.
/// </summary>
public class SkeletonModule : ModuleCore
{
	public new static string ModuleType => "SkeletonModule";
	public override string Type => ModuleType;

	public new class Commands : ModuleCore.Commands
	{
		protected Commands ( ) { }
		public const string setBones      = "SET_BONES";
		public const string setTransforms = "SET_TRANSFORMS";
	}

	private readonly List<string> _boneOrder = new ( );
	private readonly HashSet<string> _bones = new ( );
	private readonly Dictionary<string, string?> _parents = new ( );
	private readonly Dictionary<string, (double[] t, double[] r, double[] s)> _transforms = new ( );

	public BoneData[] Bones => _boneOrder
		.Select( uuid => new BoneData( uuid, _parents[ uuid ] ) )
		.ToArray( );

	public BoneTransformData[] Transforms => BoneTransforms( null );

	public SkeletonModule ( ) : this( Guid.NewGuid( ), null ) { }

	public SkeletonModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setBones, OnSetBones );
		SetOnCommand( Commands.setTransforms, OnSetTransforms );
	}

	public BoneTransformData[] BoneTransforms ( IEnumerable<string>? boneUUIDs = null )
	{
		var targets = boneUUIDs ?? _boneOrder;
		var result = new List<BoneTransformData>( );

		foreach ( var uuid in targets )
		{
			if ( !_transforms.TryGetValue( uuid, out var tr ) )
				continue;

			result.Add( new BoneTransformData(
				uuid,
				new TransformData( tr.t.ToArray( ), tr.r.ToArray( ), tr.s.ToArray( ) )
			) );
		}

		return result.ToArray( );
	}

	private static BoneData[] ParseBones ( IPayload data )
	{
		var list = new List<BoneData>( );
		foreach ( var item in data.GetArray( "bones" ) )
		{
			if ( item == null || !item.HasProperty( "UUID" ) || item.IsNull( "UUID" ) )
				continue;

			string uuid = item.GetString( "UUID" )!;
			string? parent = item.HasProperty( "parent" ) && !item.IsNull( "parent" )
				? item.GetString( "parent" )
				: null;

			list.Add( new BoneData( uuid, parent ) );
		}
		return list.ToArray( );
	}

	private static BoneTransformData[] ParseBoneTransforms ( IPayload data )
	{
		var list = new List<BoneTransformData>( );
		foreach ( var item in data.GetArray( "boneTransforms" ) )
		{
			if ( item == null || !item.HasProperty( "UUID" ) || item.IsNull( "UUID" ) ||
			     !item.HasProperty( "transform" ) || item.IsNull( "transform" ) )
				continue;

			string uuid = item.GetString( "UUID" )!;
			var tr = item.GetPayload( "transform" );
			double[]? t = tr.HasProperty( "translation" ) && !tr.IsNull( "translation" ) ? tr.GetDoubleArray( "translation" ) : null;
			double[]? r = tr.HasProperty( "rotation" ) && !tr.IsNull( "rotation" ) ? tr.GetDoubleArray( "rotation" ) : null;
			double[]? s = tr.HasProperty( "scale" ) && !tr.IsNull( "scale" ) ? tr.GetDoubleArray( "scale" ) : null;

			list.Add( new BoneTransformData( uuid, new TransformData( t, r, s ) ) );
		}
		return list.ToArray( );
	}

	private void OnSetBones ( IPayload data )
	{
		if ( data.HasProperty( "bones" ) && !data.IsNull( "bones" ) )
			SetBones( ParseBones( data ) );
	}

	private void OnSetTransforms ( IPayload data )
	{
		if ( data.HasProperty( "boneTransforms" ) && !data.IsNull( "boneTransforms" ) )
			SetTransforms( ParseBoneTransforms( data ) );
	}

	public void SetBones ( BoneData[] bones, bool sync = false )
	{
		foreach ( var bone in bones )
		{
			if ( _bones.Add( bone.UUID ) )
				_boneOrder.Add( bone.UUID );

			_parents[ bone.UUID ] = bone.parent;
			_transforms[ bone.UUID ] = (
				new double[] { 0, 0, 0 },
				new double[] { 0, 0, 0, 1 },
				new double[] { 1, 1, 1 }
			);
		}

		var allBones = Bones;
		OnChange( Commands.setBones, new { bones = allBones } );

		if ( sync )
			Output( Commands.setBones, new { bones = allBones } );
	}

	public void SetTransforms ( BoneTransformData[] boneTransforms, bool sync = false )
	{
		var updatedUUIDs = new List<string>( );

		foreach ( var entry in boneTransforms )
		{
			if ( !_transforms.TryGetValue( entry.UUID, out var tr ) )
				continue;

			updatedUUIDs.Add( entry.UUID );

			if ( entry.transform.translation != null )
			{
				for ( int i = 0; i < 3; i++ )
					tr.t[ i ] = i < entry.transform.translation.Length ? entry.transform.translation[ i ] : 0;
			}
			if ( entry.transform.rotation != null )
			{
				for ( int i = 0; i < 4; i++ )
					tr.r[ i ] = i < entry.transform.rotation.Length ? entry.transform.rotation[ i ] : 0;
			}
			if ( entry.transform.scale != null )
			{
				for ( int i = 0; i < 3; i++ )
					tr.s[ i ] = i < entry.transform.scale.Length ? entry.transform.scale[ i ] : 1;
			}
		}

		var updated = BoneTransforms( updatedUUIDs );
		OnChange( Commands.setTransforms, new { boneTransforms = updated } );

		if ( sync )
			Output( Commands.setTransforms, new { boneTransforms = updated } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "bones" ]          = Bones;
		state[ "boneTransforms" ] = Transforms;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "bones" ) && !state.IsNull( "bones" ) )
			SetBones( ParseBones( state ) );
		if ( state.HasProperty( "boneTransforms" ) && !state.IsNull( "boneTransforms" ) )
			SetTransforms( ParseBoneTransforms( state ) );
	}
}
