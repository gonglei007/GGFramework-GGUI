using System;
using System.Collections.Generic;
using UnityEngine;

namespace GGFramework.GGUI
{
    public interface IUIPrefabSource
    {
        UIPrefabLease Acquire(string name);
        IDisposable WhenAvailable(string name, Action<UIPrefabLease> ready);
        GameObject FindEffect(string name);
    }

    /// <summary>Owns a prefab and its component templates for the lifetime of an instantiated view.</summary>
    public sealed class UIPrefabLease : IDisposable
    {
        private Action release;
        public GameObject Prefab { get; }
        public IReadOnlyList<KeyValuePair<string, UIComponent>> Components { get; }

        public UIPrefabLease(GameObject prefab, Action release = null,
            IReadOnlyList<KeyValuePair<string, UIComponent>> components = null)
        {
            Prefab = prefab ? prefab : throw new ArgumentNullException(nameof(prefab));
            this.release = release;
            Components = components ?? Array.Empty<KeyValuePair<string, UIComponent>>();
        }

        public void Dispose()
        {
            var action = release;
            release = null;
            action?.Invoke();
        }
    }

    // Retains the original project's borrowed-asset behavior. Other hosts can provide owned leases.
    internal sealed class LegacyUIPrefabSource : IUIPrefabSource
    {
        public UIPrefabLease Acquire(string name)
        {
            var resources = ResourceSystem.Instance;
            return MakeLease(resources, resources.GetObject(ResourceSystem.Tag.UI, name));
        }

        public IDisposable WhenAvailable(string name, Action<UIPrefabLease> ready)
        {
            var resources = ResourceSystem.Instance;
            var lease = MakeLease(resources, resources.GetObject(ResourceSystem.Tag.UI, name));
            if (lease != null)
            {
                ready(lease);
                return null;
            }
            var group = resources.Group;
            void OnPublished(string publishedName, ResourceObject entry)
            {
                if (publishedName != name || resources.Group != group ||
                    !ReferenceEquals(resources.GetObject(ResourceSystem.Tag.UI, name), entry)) return;
                resources.ObjectPublished -= OnPublished;
                ready(MakeLease(resources, entry));
            }
            resources.ObjectPublished += OnPublished;
            return new Subscription(() => resources.ObjectPublished -= OnPublished);
        }

        public GameObject FindEffect(string name) =>
            ResourceSystem.Instance.GetObject(ResourceSystem.Tag.UI, name)?.assetObject as GameObject;

        internal static void PreloadFramework(Action<Exception> completed)
        {
            var resources = ResourceSystem.Instance;
            resources.Reset();
            resources.AddResourceItem(new ResourceItem(null, ResourceSystem.Tag.UI, "uiframework", 0));
            resources.StartLoading(completed, null);
        }

        internal static void Prioritize(string name) => ResourceSystem.Instance.ReorderDownloadListByAssetName(name);

        private static UIPrefabLease MakeLease(ResourceSystem resources, ResourceObject entry)
        {
            if (!(entry?.assetObject is GameObject prefab) || !prefab) return null;
            var templates = new List<KeyValuePair<string, UIComponent>>();
            if (prefab.GetComponent<UIPage>())
            {
                var components = resources.GetAssets<UIComponent>(ResourceSystem.Tag.UI, entry.bundleName);
                if (components != null)
                    foreach (var component in components)
                        templates.Add(new KeyValuePair<string, UIComponent>(component.assetName, component.assetObject as UIComponent));
            }
            return new UIPrefabLease(prefab, components: templates);
        }

        private sealed class Subscription : IDisposable
        {
            private Action detach;
            internal Subscription(Action detach) => this.detach = detach;
            public void Dispose()
            {
                var action = detach;
                detach = null;
                action?.Invoke();
            }
        }
    }
}
