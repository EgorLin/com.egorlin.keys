using System.Collections.Generic;
using EgorLin.Keys.Owners;
using UnityEngine;

namespace EgorLin.Keys.Collections.Data.Assets
{
	[ExecuteAlways]
	public abstract class KeyCollectionComponentBase : MonoBehaviour, IKeyCollectionContainer
	{
		public abstract IEnumerable<IKeyCollectionOwner> GetCollections();

#if UNITY_EDITOR
		private void OnEnable()
		{
			if (Application.isPlaying)
			{
				return;
			}

			foreach (var collection in GetCollections())
			{
				collection.ValidateKeys();

				if (!collection.HasOwner())
				{
					collection.SetOwner(this);
				}
			}
		}
#endif
	}
}
