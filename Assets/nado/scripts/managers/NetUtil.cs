using Unity.Netcode;

public static class NetUtil
{
    public static bool IsOffline
    {
        get
        {
            NetworkManager nm = NetworkManager.Singleton;
            return nm == null || !nm.IsListening;
        }
    }

    public static bool IsServerOrOffline
    {
        get
        {
            NetworkManager nm = NetworkManager.Singleton;
            return nm == null || !nm.IsListening || nm.IsServer;
        }
    }

    /// 
    /// Возвращает true, если это наша локальная сущность в сети (IsOwner) 
    /// ЛИБО если мы вообще играем в одиночном режиме (NetworkManager выключен).
    /// 
    public static bool IsOwnerOrOffline(NetworkBehaviour script)
    {
        if (IsOffline) return true;
        if (script == null) return false;
        return script.IsOwner;
    }

    /// 
    /// Возвращает true, если мы сервер в сети ЛИБО играем в одиночном режиме.
    /// 
    public static bool IsServerOrOfflineObj()
    {
        if (IsOffline) return true;
        NetworkManager nm = NetworkManager.Singleton;
        return nm != null && nm.IsServer;
    }
}