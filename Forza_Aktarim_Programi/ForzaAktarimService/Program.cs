using System;
using System.ServiceProcess;

namespace ForzaAktarimService
{
    static class Program
    {
        static void Main()
        {
            ServiceBase[] ServicesToRun = new ServiceBase[]
            {
                new AktarimWindowsService()
            };
            ServiceBase.Run(ServicesToRun);
        }
    }
}
