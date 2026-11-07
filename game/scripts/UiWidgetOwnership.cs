using System;
using System.Collections.Generic;

// UI rect parenting controls layout, not entity lifetime. Owners release every
// widget explicitly, in reverse creation order, before releasing their canvas.
public sealed class UiWidgetOwnership<TWidget>
{
	private readonly List<TWidget> widgets=new();
	public TWidget Own(TWidget widget) {widgets.Add(widget);return widget;}
	public void DestroyAll(Action<TWidget> destroy)
	{
		for(int i=widgets.Count-1;i>=0;i--) destroy(widgets[i]);
		widgets.Clear();
	}
}
