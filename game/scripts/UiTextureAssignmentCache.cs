using System;
using System.Collections.Generic;

// UI texture setters release/acquire native references. Keep unchanged assignments
// alive, including hidden slots, so an idle icon never reloads its image.
public sealed class UiTextureAssignmentCache<TKey> where TKey : notnull
{
	private readonly Dictionary<TKey,string> assigned=new();
	public void Assign(TKey entity,string path,Action<TKey,string> setter)
	{
		if(assigned.TryGetValue(entity,out string? previous) && previous==path) return;
		setter(entity,path);
		assigned[entity]=path;
	}
	public void Forget(TKey entity)=>assigned.Remove(entity);
	public void Clear()=>assigned.Clear();
}
