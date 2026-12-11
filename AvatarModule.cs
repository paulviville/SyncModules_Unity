#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class PoseData
{
	public double[] translation { get; }
	public double[] rotation    { get; }

	public PoseData ( double[] translation, double[] rotation )
	{
		this.translation = translation;
		this.rotation    = rotation;
	}
}

/// <summary>
/// Tracked user (VR headset and hands) placed in the scene graph.
/// Each role (head, left, right, chest) is a child ObjectModule assigned with SetParts.
/// </summary>
public class AvatarModule : ObjectModule
{
	public new static string ModuleType => "AvatarModule";
	public override string Type => ModuleType;

	public new class Commands : ObjectModule.Commands
	{
		protected Commands ( ) { }
		public const string setParts   = "SET_PARTS";
		public const string setTracked = "SET_TRACKED";
		public const string updatePose = "UPDATE_POSE";
	}

	public static class Roles
	{
		public const string head  = "head";
		public const string left  = "left";
		public const string right = "right";
		public const string chest = "chest";
	}

	public static readonly string[] TrackedRoles = { Roles.head, Roles.left, Roles.right };

	private readonly Dictionary<string, Guid?> _parts = new Dictionary<string, Guid?>
	{
		{ Roles.head,  null },
		{ Roles.left,  null },
		{ Roles.right, null },
		{ Roles.chest, null },
	};

	private readonly Dictionary<string, bool> _tracked = new Dictionary<string, bool>
	{
		{ Roles.head,  false },
		{ Roles.left,  false },
		{ Roles.right, false },
	};

	public Dictionary<string, Guid?> Parts => new Dictionary<string, Guid?>( _parts );
	public Dictionary<string, bool> Tracked => new Dictionary<string, bool>( _tracked );

	public AvatarModule ( ) : this( Guid.NewGuid( ), null ) { }

	public AvatarModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setParts, OnSetParts );
		SetOnCommand( Commands.setTracked, OnSetTracked );
		SetOnCommand( Commands.updatePose, OnUpdatePose );

		// A part removed or moved to another parent loses its role, on every peer
		SetOnChange( Commands.removeChildren, data =>
		{
			if ( data is ChildrenChangeData changed )
				ReleaseParts( changed.children );
		} );
	}

	public ObjectModule? GetPart ( string role )
	{
		if ( !_parts.TryGetValue( role, out var partUUID ) || !partUUID.HasValue )
			return null;

		return Registry?.GetModule( partUUID.Value ) as ObjectModule;
	}

	private void OnSetParts ( IPayload data )
	{
		if ( !data.HasProperty( "parts" ) || data.IsNull( "parts" ) )
			return;

		var partsPayload = data.GetPayload( "parts" );
		var parts = new Dictionary<string, Guid?>( );
		foreach ( var role in partsPayload.GetKeys( ) )
		{
			if ( partsPayload.IsNull( role ) )
			{
				parts[ role ] = null;
			}
			else
			{
				parts[ role ] = partsPayload.GetGuid( role );
			}
		}

		SetParts( parts );
	}

	private void OnSetTracked ( IPayload data )
	{
		if ( !data.HasProperty( "tracked" ) || data.IsNull( "tracked" ) )
			return;

		var trackedPayload = data.GetPayload( "tracked" );
		var tracked = new Dictionary<string, bool>( );
		foreach ( var role in trackedPayload.GetKeys( ) )
		{
			if ( !trackedPayload.IsNull( role ) )
				tracked[ role ] = trackedPayload.GetBool( role );
		}

		SetTracked( tracked );
	}

	private void OnUpdatePose ( IPayload data )
	{
		if ( !data.HasProperty( "pose" ) || data.IsNull( "pose" ) )
			return;

		var posePayload = data.GetPayload( "pose" );
		var pose = new Dictionary<string, PoseData?>( );

		foreach ( var role in TrackedRoles )
		{
			if ( !posePayload.HasProperty( role ) )
				continue;

			if ( posePayload.IsNull( role ) )
			{
				pose[ role ] = null;
			}
			else
			{
				var rolePayload = posePayload.GetPayload( role );
				double[] translation = rolePayload.GetDoubleArray( "translation" ) ?? new double[] { 0, 0, 0 };
				double[] rotation    = rolePayload.GetDoubleArray( "rotation" ) ?? new double[] { 0, 0, 0, 1 };
				pose[ role ] = new PoseData( translation, rotation );
			}
		}

		UpdatePose( pose );
	}

	public void SetParts ( Dictionary<string, Guid?> parts, bool sync = false )
	{
		var changed = new Dictionary<string, Guid?>( );

		foreach ( var kvp in parts )
		{
			string role = kvp.Key;
			Guid? partUUID = kvp.Value;

			if ( !_parts.ContainsKey( role ) )
			{
				Console.Error.WriteLine( $"AvatarModule.SetParts - unknown role {role}" );
				continue;
			}

			if ( partUUID.HasValue && !Children.Contains( partUUID.Value ) )
				AddChildren( new[] { partUUID.Value } );

			_parts[ role ] = partUUID;
			changed[ role ] = partUUID;
		}

		OnChange( Commands.setParts, new { parts = changed } );

		if ( sync )
			Output( Commands.setParts, new { parts = changed } );
	}

	public void SetTracked ( Dictionary<string, bool> tracked, bool sync = false )
	{
		var changed = new Dictionary<string, bool>( );

		foreach ( var kvp in tracked )
		{
			string role = kvp.Key;
			if ( !_tracked.ContainsKey( role ) )
				continue;

			_tracked[ role ] = kvp.Value;
			changed[ role ]  = kvp.Value;
		}

		OnChange( Commands.setTracked, new { tracked = changed } );

		if ( sync )
			Output( Commands.setTracked, new { tracked = changed } );
	}

	public void UpdatePose ( Dictionary<string, PoseData?> pose, bool sync = false )
	{
		var applied = new Dictionary<string, PoseData?>( );
		var tracked = new Dictionary<string, bool>( );

		foreach ( var role in TrackedRoles )
		{
			if ( !pose.TryGetValue( role, out var rolePose ) )
				continue;

			if ( rolePose == null )
			{
				applied[ role ] = null;
				tracked[ role ] = false;
				continue;
			}

			var poseCopy = new PoseData( rolePose.translation.ToArray( ), rolePose.rotation.ToArray( ) );
			applied[ role ] = poseCopy;
			tracked[ role ] = true;

			GetPart( role )?.UpdateTransform( new TransformData( poseCopy.translation, poseCopy.rotation ) );
		}

		if ( applied.TryGetValue( Roles.head, out var headPose ) && headPose != null )
		{
			var chestPose = ChestPose( headPose );
			GetPart( Roles.chest )?.UpdateTransform( new TransformData( chestPose.translation, chestPose.rotation ) );
		}

		bool trackedChanged = tracked.Any( kvp => kvp.Value != _tracked[ kvp.Key ] );
		if ( trackedChanged )
			SetTracked( tracked );

		OnChange( Commands.updatePose, new { pose = applied } );

		if ( sync )
			Output( Commands.updatePose, new { pose = applied } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "parts" ]   = Parts;
		state[ "tracked" ] = Tracked;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "parts" ) && !state.IsNull( "parts" ) )
			OnSetParts( state );
		if ( state.HasProperty( "tracked" ) && !state.IsNull( "tracked" ) )
			OnSetTracked( state );
	}

	public static PoseData ChestPose ( PoseData head )
	{
		double x = head.rotation[ 0 ];
		double y = head.rotation[ 1 ];
		double z = head.rotation[ 2 ];
		double w = head.rotation[ 3 ];

		double backX = 2.0 * ( x * z + w * y );
		double backZ = 1.0 - 2.0 * ( x * x + y * y );
		double yaw = Math.Atan2( backX, backZ );

		return new PoseData(
			head.translation.ToArray( ),
			new double[] { 0, Math.Sin( yaw / 2.0 ), 0, Math.Cos( yaw / 2.0 ) }
		);
	}

	private void ReleaseParts ( Guid[] removedChildren )
	{
		var released = new Dictionary<string, Guid?>( );
		foreach ( var kvp in _parts )
		{
			if ( kvp.Value.HasValue && removedChildren.Contains( kvp.Value.Value ) )
				released[ kvp.Key ] = null;
		}

		if ( released.Count > 0 )
			SetParts( released );
	}
}
