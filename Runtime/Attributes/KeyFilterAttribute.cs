using System;
using UnityEngine;

namespace EgorLin.Keys.Attributes
{
	[AttributeUsage(AttributeTargets.Field, AllowMultiple = false, Inherited = true)]
	public sealed class KeyFilterAttribute : PropertyAttribute
	{
		public string PathPrefix { get; }
		public Type ContainerType { get; }

		public KeyFilterAttribute(string pathPrefix)
		{
			PathPrefix = pathPrefix ?? string.Empty;
		}

		public KeyFilterAttribute(Type containerType)
		{
			ContainerType = containerType;
		}
	}
}
