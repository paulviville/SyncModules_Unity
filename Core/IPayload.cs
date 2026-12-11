#nullable enable
using System;

public interface IPayload
{
	string?     GetString           ( string property );
	double      GetDouble           ( string property );
	bool        GetBool             ( string property );
	double[]?   GetDoubleArray      ( string property );
	double[][]? GetDoubleArrayArray ( string property );
	string[]?   GetStringArray      ( string property );
	Guid        GetGuid             ( string property );
	bool        HasProperty         ( string property );
	bool        IsNull              ( string property );
	string[]    GetKeys             ( );
	IPayload    GetPayload          ( string property );
	IPayload?[] GetArray            ( string property );
	object?     GetValue            ( string property );
}
