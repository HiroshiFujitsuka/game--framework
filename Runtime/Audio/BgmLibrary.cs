using System.Collections.Generic;

namespace GameBase.Audio
{
    /// <summary>
    /// 登録されたBGMカタログをまとめて検索するライブラリ。
    /// 同じカタログを複数回登録でき、登録した回数だけ解除するまで残る。
    /// </summary>
    public sealed class BgmLibrary
    {
        private readonly List<Registration> _registrations = new List<Registration>();

        internal void Add(BgmCatalog catalog, object owner)
        {
            if (catalog != null)
            {
                _registrations.Add(new Registration(catalog, owner));
            }
        }

        internal void Remove(BgmCatalog catalog, object owner)
        {
            for (var i = _registrations.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(_registrations[i].Owner, owner) && _registrations[i].Catalog == catalog)
                {
                    _registrations.RemoveAt(i);
                    return;
                }
            }
        }

        /// <summary>
        /// 後から登録されたカタログを優先して、指定したIDのエントリーを探す。
        /// </summary>
        /// <param name="id">BGMのID。</param>
        /// <returns>見つかったエントリー。見つからない場合は null。</returns>
        public BgmCatalog.Entry Find(string id)
        {
            for (var i = _registrations.Count - 1; i >= 0; i--)
            {
                BgmCatalog.Entry entry = _registrations[i].Catalog.Find(id);
                if (entry != null)
                {
                    return entry;
                }
            }

            return null;
        }

        private readonly struct Registration
        {
            public Registration(BgmCatalog catalog, object owner)
            {
                Catalog = catalog;
                Owner = owner;
            }

            public BgmCatalog Catalog { get; }

            public object Owner { get; }
        }
    }
}
