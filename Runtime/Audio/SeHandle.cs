namespace GameBase.Audio
{
    /// <summary>
    /// 再生中のSEを指すハンドル。チャンネル番号と世代番号で、再利用された別のSEを止めないようにする。
    /// default のハンドルは何も指さない。
    /// </summary>
    public readonly struct SeHandle
    {
        internal SeHandle(int channel, int version)
        {
            Channel = channel;
            Version = version;
        }

        internal int Channel { get; }

        internal int Version { get; }
    }
}
