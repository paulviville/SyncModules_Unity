#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class ChildrenChangeData
{
	public Guid[] children { get; }

	public ChildrenChangeData ( Guid[] children )
	{
		this.children = children;
	}
}

/// <summary>
/// Node of the scene graph: a transform with a parent and children.
/// Children are other ObjectModules of the same registry, by UUID.
/// A module without parent has the root UUID (Guid.Empty) as parent.
/// </summary>
public class ObjectModule : TransformModule
{
	public static readonly Guid RootUUID = Guid.Empty;

	public new static string ModuleType => "ObjectModule";
	public override string Type => ModuleType;

	public new class Commands : TransformModule.Commands
	{
		protected Commands ( ) { }
		public const string addChildren    = "ADD_CHILDREN";
		public const string removeChildren = "REMOVE_CHILDREN";
	}

	/// <summary>
	/// Local changes, not commands: notified with SetOnChange, never sent.
	/// </summary>
	public class Changes
	{
		protected Changes ( ) { }
		public const string setParent = "SET_PARENT";
	}

	private Guid _parent = RootUUID;
	private readonly List<Guid> _children = new ( );
	private readonly HashSet<Guid> _childrenSet = new ( );

	public Guid Parent => _parent;
	public Guid[] Children => _children.ToArray( );
	public bool IsObject => true;

	public ObjectModule ( ) : this( Guid.NewGuid( ), null ) { }

	public ObjectModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.addChildren, OnAddChildren );
		SetOnCommand( Commands.removeChildren, OnRemoveChildren );
	}

	internal void SetParentInternal ( Guid parentUUID )
	{
		if ( parentUUID == _parent )
			return;

		_parent = parentUUID;
		OnChange( Changes.setParent, new { parent = parentUUID } );
	}

	private void OnAddChildren ( IPayload data )
	{
		if ( !data.HasProperty( "children" ) || data.IsNull( "children" ) )
			return;

		string[]? raw = data.GetStringArray( "children" );
		if ( raw == null )
			return;

		var parsed = new List<Guid>( );
		foreach ( var s in raw )
		{
			if ( Guid.TryParse( s, out var guid ) )
				parsed.Add( guid );
		}

		AddChildren( parsed );
	}

	private void OnRemoveChildren ( IPayload data )
	{
		if ( !data.HasProperty( "children" ) || data.IsNull( "children" ) )
			return;

		string[]? raw = data.GetStringArray( "children" );
		if ( raw == null )
			return;

		var parsed = new List<Guid>( );
		foreach ( var s in raw )
		{
			if ( Guid.TryParse( s, out var guid ) )
				parsed.Add( guid );
		}

		RemoveChildren( parsed );
	}

	public void AddChildren ( IEnumerable<Guid> children, bool sync = false )
	{
		var addedChildren = new List<Guid>( );

		foreach ( var child in children )
		{
			if ( child == UUID || IsAncestor( child ) )
				continue;

			if ( !( Registry?.GetModule( child ) is ObjectModule module ) )
				continue;

			if ( module.Parent != RootUUID && module.Parent != UUID )
			{
				if ( Registry?.GetModule( module.Parent ) is ObjectModule previousParent )
					previousParent.DetachChild( child );
			}

			module.SetParentInternal( UUID );
			addedChildren.Add( child );
			if ( _childrenSet.Add( child ) )
				_children.Add( child );
		}

		var addedArray = addedChildren.ToArray( );
		var changeData = new ChildrenChangeData( addedArray );
		OnChange( Commands.addChildren, changeData );

		if ( sync )
			Output( Commands.addChildren, changeData );
	}

	public void RemoveChildren ( IEnumerable<Guid> children, bool sync = false )
	{
		var removedChildren = new List<Guid>( );

		foreach ( var child in children )
		{
			if ( !_childrenSet.Contains( child ) )
				continue;

			if ( Registry?.GetModule( child ) is ObjectModule module )
				module.SetParentInternal( RootUUID );

			removedChildren.Add( child );
			_childrenSet.Remove( child );
			_children.Remove( child );
		}

		var removedArray = removedChildren.ToArray( );
		var changeData = new ChildrenChangeData( removedArray );
		OnChange( Commands.removeChildren, changeData );

		if ( sync )
			Output( Commands.removeChildren, changeData );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "children" ] = Children;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "children" ) && !state.IsNull( "children" ) )
			OnAddChildren( state );
	}

	public override void Delete ( bool sync = false )
	{
		if ( Parent != RootUUID )
		{
			if ( Registry?.GetModule( Parent ) is ObjectModule parentModule )
				parentModule.RemoveChildren( new[] { UUID }, sync );
		}

		RemoveChildren( Children, sync );

		base.Delete( sync );
	}

	private void DetachChild ( Guid child )
	{
		if ( _childrenSet.Remove( child ) )
		{
			_children.Remove( child );
			OnChange( Commands.removeChildren, new ChildrenChangeData( new[] { child } ) );
		}
	}

	private bool IsAncestor ( Guid targetUUID )
	{
		var visited = new HashSet<Guid>( );
		Guid current = _parent;
		while ( current != RootUUID && !visited.Contains( current ) )
		{
			if ( current == targetUUID )
				return true;

			visited.Add( current );
			if ( Registry?.GetModule( current ) is ObjectModule currentModule )
				current = currentModule.Parent;
			else
				break;
		}
		return false;
	}
}
