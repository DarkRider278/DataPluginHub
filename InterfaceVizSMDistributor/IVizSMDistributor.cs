namespace InterfaceVizSMDistributor
{
    public interface IVizSMDistributor
    {
        bool SendData(int pool, string key, string value);
    }
}
