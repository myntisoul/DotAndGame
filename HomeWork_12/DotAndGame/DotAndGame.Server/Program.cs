using DotAndGame.Server;

var server = new TcpGameServer();
await server.RunAsync(8888);
