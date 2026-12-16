#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

public class NodeMapEntry
{
	public int    nodeId   { get; }
	public string nodeUUID { get; }

	public NodeMapEntry ( int nodeId, string nodeUUID )
	{
		this.nodeId   = nodeId;
		this.nodeUUID = nodeUUID;
	}

	public NodeMapEntry ( int nodeId, Guid nodeUUID )
		: this( nodeId, nodeUUID.ToString( ) ) { }
}

public class SceneGraphNodeData
{
	public string         UUID      { get; }
	public string?        parent    { get; }
	public string[]?      children  { get; }
	public TransformData? transform { get; }
	public bool?          locked    { get; }

	public SceneGraphNodeData (
		string UUID,
		string? parent = null,
		string[]? children = null,
		TransformData? transform = null,
		bool? locked = null )
	{
		this.UUID      = UUID;
		this.parent    = parent;
		this.children  = children;
		this.transform = transform;
		this.locked    = locked;
	}
}

/// <summary>
/// Node hierarchy, transforms and lock flags of a GLTFModule, not synchronized by itself.
/// Legacy, kept for compatibility.
/// </summary>
public class SceneGraph
{
	public const string RootUUID = "00000000-0000-0000-0000-000000000000";

	private readonly List<string> _nodeOrder = new ( );
	private readonly HashSet<string> _nodes = new ( );
	private readonly HashSet<string> _roots = new ( );
	private readonly Dictionary<string, string> _parent = new ( );
	private readonly Dictionary<string, List<string>> _children = new ( );
	private readonly Dictionary<string, (double[] t, double[] r, double[] s)> _transform = new ( );
	private readonly Dictionary<string, bool> _locked = new ( );

	public string[] NodeUUIDs => _nodeOrder.ToArray( );
	public SceneGraphNodeData[] Nodes => NodesData( _nodeOrder );

	public void AddNode ( SceneGraphNodeData node )
	{
		string uuid = node.UUID;
		if ( _nodes.Add( uuid ) )
			_nodeOrder.Add( uuid );

		if ( !_parent.ContainsKey( uuid ) )
		{
			_parent[ uuid ] = node.parent ?? RootUUID;
			_roots.Add( uuid );
		}

		var childList = new List<string>( );
		if ( node.children != null )
		{
			foreach ( var childUUID in node.children )
			{
				if ( !childList.Contains( childUUID ) )
					childList.Add( childUUID );
				_parent[ childUUID ] = uuid;
				_roots.Remove( childUUID );
			}
		}
		_children[ uuid ] = childList;

		var t = new double[] { 0, 0, 0 };
		var r = new double[] { 0, 0, 0, 1 };
		var s = new double[] { 1, 1, 1 };

		if ( node.transform?.translation != null )
		{
			for ( int i = 0; i < 3; i++ )
				t[ i ] = i < node.transform.translation.Length ? node.transform.translation[ i ] : 0;
		}
		if ( node.transform?.rotation != null )
		{
			for ( int i = 0; i < 4; i++ )
				r[ i ] = i < node.transform.rotation.Length ? node.transform.rotation[ i ] : 0;
		}
		if ( node.transform?.scale != null )
		{
			for ( int i = 0; i < 3; i++ )
				s[ i ] = i < node.transform.scale.Length ? node.transform.scale[ i ] : 1;
		}

		_transform[ uuid ] = ( t, r, s );
		_locked[ uuid ] = node.locked ?? false;
	}

	public void UpdateNode ( SceneGraphNodeData node )
	{
		string uuid = node.UUID;
		if ( !_nodes.Contains( uuid ) )
			return;

		if ( !string.IsNullOrEmpty( node.parent ) )
			_parent[ uuid ] = node.parent!;

		if ( node.children != null )
			_children[ uuid ] = node.children.Distinct( ).ToList( );

		if ( node.transform != null && _transform.TryGetValue( uuid, out var existing ) )
		{
			if ( node.transform.translation != null )
			{
				for ( int i = 0; i < 3; i++ )
					existing.t[ i ] = i < node.transform.translation.Length ? node.transform.translation[ i ] : 0;
			}
			if ( node.transform.rotation != null )
			{
				for ( int i = 0; i < 4; i++ )
					existing.r[ i ] = i < node.transform.rotation.Length ? node.transform.rotation[ i ] : 0;
			}
			if ( node.transform.scale != null )
			{
				for ( int i = 0; i < 3; i++ )
					existing.s[ i ] = i < node.transform.scale.Length ? node.transform.scale[ i ] : 1;
			}
		}

		if ( node.locked.HasValue )
			_locked[ uuid ] = node.locked.Value;
	}

	public TransformData? NodeTransform ( string nodeUUID )
	{
		if ( !_transform.TryGetValue( nodeUUID, out var tr ) )
			return null;

		return new TransformData( tr.t.ToArray( ), tr.r.ToArray( ), tr.s.ToArray( ) );
	}

	public string? NodeParent ( string nodeUUID )
	{
		return _parent.TryGetValue( nodeUUID, out var p ) ? p : null;
	}

	public string[] NodeChildren ( string nodeUUID )
	{
		return _children.TryGetValue( nodeUUID, out var c ) ? c.ToArray( ) : Array.Empty<string>( );
	}

	public bool NodeLocked ( string nodeUUID )
	{
		return _locked.TryGetValue( nodeUUID, out var l ) && l;
	}

	public SceneGraphNodeData[] NodesData ( IEnumerable<string> nodeUUIDs )
	{
		var nodes = new List<SceneGraphNodeData>( );
		foreach ( var uuid in nodeUUIDs )
		{
			if ( !_nodes.Contains( uuid ) )
				continue;

			nodes.Add( new SceneGraphNodeData(
				uuid,
				NodeParent( uuid ),
				NodeChildren( uuid ),
				NodeTransform( uuid ),
				NodeLocked( uuid )
			) );
		}
		return nodes.ToArray( );
	}

	public void Clear ( )
	{
		_nodeOrder.Clear( );
		_nodes.Clear( );
		_roots.Clear( );
		_parent.Clear( );
		_children.Clear( );
		_transform.Clear( );
		_locked.Clear( );
	}

	public void LockNode ( string nodeUUID ) => _locked[ nodeUUID ] = true;
	public void UnlockNode ( string nodeUUID ) => _locked[ nodeUUID ] = false;

	public bool Locked ( string nodeUUID )
	{
		bool isLocked = NodeLocked( nodeUUID );

		var visited = new HashSet<string>( );
		string? parentUUID = NodeParent( nodeUUID );
		while ( parentUUID != null && parentUUID != RootUUID && visited.Add( parentUUID ) )
		{
			isLocked |= NodeLocked( parentUUID );
			parentUUID = NodeParent( parentUUID );
		}

		var queue = new Queue<string>( NodeChildren( nodeUUID ) );
		var visitedChildren = new HashSet<string>( );
		while ( queue.Count > 0 )
		{
			string childUUID = queue.Dequeue( );
			if ( !visitedChildren.Add( childUUID ) )
				continue;
			isLocked |= NodeLocked( childUUID );
			foreach ( var grandChild in NodeChildren( childUUID ) )
				queue.Enqueue( grandChild );
		}

		return isLocked;
	}
}

/// <summary>
/// glTF file with synchronized node transforms and a lock.
/// Legacy, kept for compatibility.
/// </summary>
public class GLTFModule : FileModule
{
	public const string RootUUID = SceneGraph.RootUUID;

	public new static string ModuleType => "GLTFModule";
	public override string Type => ModuleType;

	public new class Commands : FileModule.Commands
	{
		protected Commands ( ) { }
		public const string setSceneGraph = "SET_SCENE_GRAPH";
		public const string setNodes      = "SET_NODES";
		public const string updateNodes   = "UPDATE_NODES";
		public const string setNodesMap   = "SET_NODES_MAP";
		public const string clear         = "CLEAR";
		public const string @lock         = "LOCK";
	}

	private readonly SceneGraph _sceneGraph = new ( );
	private readonly Dictionary<int, string> _nodesMap = new ( );
	private readonly List<int> _nodesMapOrder = new ( );

	public string[] NodeUUIDs => _sceneGraph.NodeUUIDs;
	public SceneGraphNodeData[] Nodes => _sceneGraph.Nodes;
	public NodeMapEntry[] NodesMap => _nodesMapOrder.Select( id => new NodeMapEntry( id, _nodesMap[ id ] ) ).ToArray( );

	public GLTFModule ( ) : this( Guid.NewGuid( ), null ) { }

	public GLTFModule ( Guid UUID, string? label = null ) : base( UUID, label )
	{
		SetOnCommand( Commands.setNodes, OnSetNodes );
		SetOnCommand( Commands.updateNodes, OnUpdateNodes );
		SetOnCommand( Commands.setNodesMap, OnSetNodesMap );
		SetOnCommand( Commands.@lock, OnLock );
	}

	public TransformData? NodeTransform ( string nodeUUID ) => _sceneGraph.NodeTransform( nodeUUID );

	private static SceneGraphNodeData[] ParseNodes ( IPayload data )
	{
		var result = new List<SceneGraphNodeData>( );
		foreach ( var item in data.GetArray( "nodes" ) )
		{
			if ( item == null || !item.HasProperty( "UUID" ) || item.IsNull( "UUID" ) )
				continue;

			string uuid = item.GetString( "UUID" )!;
			string? parent = item.HasProperty( "parent" ) && !item.IsNull( "parent" )
				? item.GetString( "parent" )
				: null;
			string[]? children = item.HasProperty( "children" ) && !item.IsNull( "children" )
				? item.GetStringArray( "children" )
				: null;

			TransformData? transform = null;
			if ( item.HasProperty( "transform" ) && !item.IsNull( "transform" ) )
			{
				var tPayload = item.GetPayload( "transform" );
				double[]? t = tPayload.HasProperty( "translation" ) && !tPayload.IsNull( "translation" ) ? tPayload.GetDoubleArray( "translation" ) : null;
				double[]? r = tPayload.HasProperty( "rotation" ) && !tPayload.IsNull( "rotation" ) ? tPayload.GetDoubleArray( "rotation" ) : null;
				double[]? s = tPayload.HasProperty( "scale" ) && !tPayload.IsNull( "scale" ) ? tPayload.GetDoubleArray( "scale" ) : null;
				transform = new TransformData( t, r, s );
			}

			bool? locked = item.HasProperty( "locked" ) && !item.IsNull( "locked" )
				? item.GetBool( "locked" )
				: (bool?)null;

			result.Add( new SceneGraphNodeData( uuid, parent, children, transform, locked ) );
		}
		return result.ToArray( );
	}

	private static NodeMapEntry[] ParseNodesMap ( IPayload data )
	{
		var result = new List<NodeMapEntry>( );
		foreach ( var item in data.GetArray( "nodesMap" ) )
		{
			if ( item == null || !item.HasProperty( "nodeId" ) || item.IsNull( "nodeId" ) ||
			     !item.HasProperty( "nodeUUID" ) || item.IsNull( "nodeUUID" ) )
				continue;

			object? rawId = item.GetValue( "nodeId" );
			int nodeId = rawId is string strId ? int.Parse( strId ) : Convert.ToInt32( rawId );
			string nodeUUID = item.GetString( "nodeUUID" )!;
			result.Add( new NodeMapEntry( nodeId, nodeUUID ) );
		}
		return result.ToArray( );
	}

	private void OnSetNodes ( IPayload data )
	{
		if ( data.HasProperty( "nodes" ) && !data.IsNull( "nodes" ) )
			SetNodes( ParseNodes( data ) );
	}

	private void OnUpdateNodes ( IPayload data )
	{
		if ( data.HasProperty( "nodes" ) && !data.IsNull( "nodes" ) )
			UpdateNodes( ParseNodes( data ) );
	}

	private void OnSetNodesMap ( IPayload data )
	{
		if ( data.HasProperty( "nodesMap" ) && !data.IsNull( "nodesMap" ) )
			SetNodesMap( ParseNodesMap( data ) );
	}

	private void OnLock ( IPayload data )
	{
		if ( data.HasProperty( "lock" ) && !data.IsNull( "lock" ) )
			SetLock( data.GetBool( "lock" ) );
	}

	public void SetNodesMap ( NodeMapEntry[] nodesMap, bool sync = false )
	{
		foreach ( var entry in nodesMap )
		{
			if ( !_nodesMap.ContainsKey( entry.nodeId ) )
				_nodesMapOrder.Add( entry.nodeId );
			_nodesMap[ entry.nodeId ] = entry.nodeUUID;
		}

		OnChange( Commands.setNodesMap, new { nodesMap } );

		if ( sync )
			Output( Commands.setNodesMap, new { nodesMap } );
	}

	public void SetNodes ( SceneGraphNodeData[] nodes, bool sync = false )
	{
		var nodeUUIDs = new List<string>( );
		foreach ( var node in nodes )
		{
			_sceneGraph.AddNode( node );
			nodeUUIDs.Add( node.UUID );
		}

		var nodesData = _sceneGraph.NodesData( nodeUUIDs );
		OnChange( Commands.setNodes, new { nodes = nodesData } );

		if ( sync )
			Output( Commands.setNodes, new { nodes = nodesData } );
	}

	public void UpdateNodes ( SceneGraphNodeData[] nodes, bool sync = false )
	{
		var nodeUUIDs = new List<string>( );
		foreach ( var node in nodes )
		{
			_sceneGraph.UpdateNode( node );
			nodeUUIDs.Add( node.UUID );
		}

		var nodesData = _sceneGraph.NodesData( nodeUUIDs );
		OnChange( Commands.updateNodes, new { nodes = nodesData } );

		if ( sync )
			Output( Commands.updateNodes, new { nodes = nodesData } );
	}

	/// <summary>
	/// Stored by ModuleCore (notifies Commands.setLock too), sent as LOCK for compatibility.
	/// </summary>
	public override void SetLock ( bool @lock, bool sync = false )
	{
		base.SetLock( @lock, false );

		OnChange( Commands.@lock, new { @lock = Lock } );

		if ( sync )
			Output( Commands.@lock, new { @lock = Lock } );
	}

	public override Dictionary<string, object?> GetState ( )
	{
		var state = base.GetState( );
		state[ "nodesMap" ] = NodesMap;
		state[ "nodes" ]    = Nodes;
		return state;
	}

	public override void SetState ( IPayload state )
	{
		base.SetState( state );
		if ( state.HasProperty( "nodesMap" ) && !state.IsNull( "nodesMap" ) )
			SetNodesMap( ParseNodesMap( state ), false );
		if ( state.HasProperty( "nodes" ) && !state.IsNull( "nodes" ) )
			SetNodes( ParseNodes( state ), false );
	}
}
