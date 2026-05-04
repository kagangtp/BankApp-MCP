namespace StandaloneMcpServer.Helpers;

public static class BannerHelper
{
    public static void PrintLogo()
    {
        var banner = """
            ____              __   ___                __  _____________ 
           / __ )____ _____  / /__/   |  ____  ____  /  |/  / ____/ __ \
          / __  / __ `/ __ \/ //_/ /| | / __ \/ __ \/ /|_/ / /   / /_/ /
         / /_/ / /_/ / / / / ,< / ___ |/ /_/ / /_/ / /  / / /___/ ____/ 
        /_____/\__,_/_/ /_/_/|_/_/  |_/ .___/ .___/_/  /_/\____/_/      
                                     /_/   /_/                          
        """;

        Console.WriteLine(banner);
    }
}
