using System.Collections.Generic;

namespace GameBase.Audio
{
    /// <summary>
    /// 登録されたBGMカタログをまとめて検索するライブラリ。
    /// 同じカタログを複数回登録でき、登録した回数だけ解除するまで残る。
    /// </summary>
    public sealed class BgmLibrary
    {
        private readonly List<BgmCatalog> _catalogs = new List<BgmCatalog>();

        internal void Add(BgmCatalog catalog)
        {
            if (catalog != null)
            {
                _catalogs.Add(catalog);
            }
        }

        internal void Remove(BgmCatalog catalog)
        {
            _catalogs.Remove(catalog);
        }

        /// <summary>
        /// 後から登録されたカタログを優先して、指定したIDのエントリーを探す。
        /// </summary>
        /// <param name="id">BGMのID。</param>
        /// <returns>見つかったエントリー。見つからない場合は null。</returns>
        public BgmCatalog.Entry Find(string id)
        {
            for (var i = _catalogs.Count - 1; i >= 0; i--)
            {
                BgmCatalog.Entry entry = _catalogs[i].Find(id);
                if (entry != null)
                {
                    return entry;
                }
            }

            return null;
        }
    }
}
