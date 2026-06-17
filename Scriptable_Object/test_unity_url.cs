using System;
using System.Net;

class Program {
    static void Main() {
        string url1 = "https://images.unsplash.com/photo-1658999185075-3d24b187643f?q=80&w=3270&auto=format&fit=crop&ixlib=rb-4.1.0&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8fGVufDB8fHx8fA==";
        string url2 = "https://images.unsplash.com/photo-1658999185075-3d24b187643f?q=80&w=3270&auto=format&fit=crop&ixlib=rb-4.1.0&ixid=M3wxMjA3fDB8MHxwaG90by1wYWdlfHx8fGVufDB8fHx8fA%3D%3D";
        
        Console.WriteLine("Original 1: " + url1);
        Console.WriteLine("Escaped 1: " + Uri.EscapeUriString(url1));
        
        Console.WriteLine("Original 2: " + url2);
        Console.WriteLine("Escaped 2: " + Uri.EscapeUriString(url2));
    }
}
