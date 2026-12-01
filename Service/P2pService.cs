using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using BlockChain1.Models;

namespace BlockChain1.Service
{
    public class P2pService
    {
        private readonly BlockChain chain;
        private readonly TcpListener listener;
        private readonly int selfPort;
        private readonly List<(string ip, int port)> connectedPeers = new List<(string ip, int port)>();
        private readonly HashSet<string> seenTransactionIds = new HashSet<string>();

        public IReadOnlyList<(string ip, int port)> Peers => connectedPeers.AsReadOnly();

        public P2pService(BlockChain chain, int port)
        {
            this.chain = chain;
            selfPort = port;
            listener = new TcpListener(IPAddress.Loopback, port);
        }

        public void AddPeer(string ip, int port)
        {
            if (string.IsNullOrWhiteSpace(ip) || port <= 0)
            {
                return;
            }

            if ((ip == "127.0.0.1" || ip == IPAddress.Loopback.ToString()) && port == selfPort)
            {
                return;
            }

            lock (connectedPeers)
            {
                if (!connectedPeers.Contains((ip, port)))
                {
                    connectedPeers.Add((ip, port));
                }
            }
        }

        private List<(string ip, int port)> GetKnownPeersSnapshot(int? requesterPort = null)
        {
            lock (connectedPeers)
            {
                var result = new List<(string ip, int port)>(connectedPeers);
                var selfPeer = ("127.0.0.1", selfPort);
                if (!result.Contains(selfPeer))
                {
                    result.Add(selfPeer);
                }

                if (requesterPort.HasValue)
                {
                    result.RemoveAll(p => p.port == requesterPort.Value &&
                        (p.ip == "127.0.0.1" || p.ip == IPAddress.Loopback.ToString()));
                }

                return result;
            }
        }

        public async Task SyncPeersAsync()
        {
            List<(string ip, int port)> targets;
            lock (connectedPeers)
            {
                targets = new List<(string ip, int port)>(connectedPeers);
            }

            foreach (var peer in targets)
            {
                try
                {
                    using var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(peer.ip, peer.port);

                    using var networkStream = tcpClient.GetStream();
                    using var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    };
                    using var reader = new StreamReader(networkStream, Encoding.UTF8, leaveOpen: true);

                    var requestMessage = new NetworkMessage
                    {
                        Type = "GET_PEERS",
                        Data = JsonSerializer.SerializeToElement(selfPort)
                    };
                    var jsonRequest = JsonSerializer.Serialize(requestMessage);
                    await writer.WriteLineAsync(jsonRequest);

                    var jsonResponse = await reader.ReadLineAsync();
                    if (jsonResponse == null)
                    {
                        continue;
                    }

                    var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(jsonResponse);
                    if (responseMessage?.Type == "PEERS")
                    {
                        var receivedPeers = responseMessage.Data.Deserialize<List<PeerInfo>>();
                        if (receivedPeers == null)
                        {
                            continue;
                        }

                        int addedCount = 0;
                        foreach (var p in receivedPeers)
                        {
                            int beforeCount;
                            lock (connectedPeers)
                            {
                                beforeCount = connectedPeers.Count;
                            }

                            AddPeer(p.Ip, p.Port);

                            lock (connectedPeers)
                            {
                                if (connectedPeers.Count > beforeCount)
                                {
                                    addedCount++;
                                }
                            }
                        }

                        if (addedCount > 0)
                        {
                            Console.WriteLine($"Discovered {addedCount} new peers {peer.ip}:{peer.port}");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while syncing peers with {peer.ip}:{peer.port}. Error: {ex.Message}");
                }
            }
        }

        public async Task BroadcastTransaction(Transaction transaction)
        {
            if (transaction == null)
            {
                return;
            }

            lock (seenTransactionIds)
            {
                seenTransactionIds.Add(transaction.Id);
            }

            var message = new NetworkMessage
            {
                Type = "TRANSACTION",
                Data = JsonSerializer.SerializeToElement(transaction)
            };
            var jsonMessage = JsonSerializer.Serialize(message);

            List<(string ip, int port)> targets;
            lock (connectedPeers)
            {
                targets = new List<(string ip, int port)>(connectedPeers);
            }

            foreach (var peer in targets)
            {
                try
                {
                    using var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(peer.ip, peer.port);

                    using var networkStream = tcpClient.GetStream();
                    using var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    };
                    await writer.WriteLineAsync(jsonMessage);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while broadcasting transaction to {peer.ip}:{peer.port}. Error: {ex.Message}");
                }
            }
        }

        public async Task BroadcastBlock(Block block)
        {
            var message = new NetworkMessage
            {
                Type = "BLOCK",
                Data = JsonSerializer.SerializeToElement(block)
            };
            var jsonMessage = JsonSerializer.Serialize(message);

            List<(string ip, int port)> targets;
            lock (connectedPeers)
            {
                targets = new List<(string ip, int port)>(connectedPeers);
            }

            foreach (var peer in targets)
            {
                try
                {
                    using var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(peer.ip, peer.port);

                    using var networkStream = tcpClient.GetStream();
                    using var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    };
                    await writer.WriteLineAsync(jsonMessage);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while broadcasting block to {peer.ip}:{peer.port}. Error: {ex.Message}");
                }
            }
        }
        public async Task BroadcastBlockByIndexAsync(int index)
        {
            Block? block;
            lock (chain)
            {
                block = chain.GetBlockByIndex(index);
            }

            if (block == null)
            {
                Console.WriteLine($"Block with index {index} was not found in local chain.");
                return;
            }

            Console.WriteLine($"Re-broadcasting block #{block.Index}...");
            await BroadcastBlock(block);
        }

        public async Task RequestBlockByIndexAsync(int index)
        {
            List<(string ip, int port)> targets;
            lock (connectedPeers)
            {
                targets = new List<(string ip, int port)>(connectedPeers);
            }

            foreach (var peer in targets)
            {
                try
                {
                    using var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(peer.ip, peer.port);

                    using var networkStream = tcpClient.GetStream();
                    using var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    };
                    using var reader = new StreamReader(networkStream, Encoding.UTF8, leaveOpen: true);

                    var requestMessage = new NetworkMessage
                    {
                        Type = "GET_BLOCK",
                        Data = JsonSerializer.SerializeToElement(index)
                    };
                    await writer.WriteLineAsync(JsonSerializer.Serialize(requestMessage));

                    var jsonResponse = await reader.ReadLineAsync();
                    if (jsonResponse == null)
                    {
                        continue;
                    }

                    var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(jsonResponse);
                    if (responseMessage?.Type == "BLOCK")
                    {
                        var receivedBlock = responseMessage.Data.Deserialize<Block>();
                        if (receivedBlock != null)
                        {
                            bool added = false;
                            lock (chain)
                            {
                                added = chain.TryAddBlock(receivedBlock);
                                if (added)
                                {
                                    chain.RegisterBlockTransactionHashes(receivedBlock);
                                }
                            }

                            if (added)
                            {
                                Console.WriteLine($"Recovered and added block #{receivedBlock.Index} from {peer.ip}:{peer.port}");
                                return;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error requesting block #{index} from {peer.ip}:{peer.port}. Error: {ex.Message}");
                }
            }
        }

        public async Task SyncChainAsync()
        {
            await SyncPeersAsync();

            List<(string ip, int port)> targets;
            lock (connectedPeers)
            {
                targets = new List<(string ip, int port)>(connectedPeers);
            }

            foreach (var peer in targets)
            {
                try
                {
                    using var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(peer.ip, peer.port);

                    using var networkStream = tcpClient.GetStream();
                    using var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    };
                    using var reader = new StreamReader(networkStream, Encoding.UTF8, leaveOpen: true);

                    var requestMessage = new NetworkMessage { Type = "GET_CHAIN" };
                    var jsonRequest = JsonSerializer.Serialize(requestMessage);
                    await writer.WriteLineAsync(jsonRequest);

                    var jsonResponse = await reader.ReadLineAsync();
                    if (jsonResponse == null)
                    {
                        continue;
                    }

                    var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(jsonResponse);
                    if (responseMessage?.Type == "CHAIN")
                    {
                        var receivedChain = responseMessage.Data.Deserialize<List<Block>>();
                        if (receivedChain == null)
                        {
                            continue;
                        }

                        bool replaced;
                        lock (chain)
                        {
                            replaced = chain.TryReplaceChain(receivedChain);
                            if (replaced)
                            {
                                foreach (var block in chain.Chain)
                                {
                                    chain.RegisterBlockTransactionHashes(block);
                                }
                            }
                        }

                        Console.WriteLine(replaced
                            ? $"Chain synchronized with peer {peer.ip}:{peer.port}"
                            : $"Local chain kept (peer {peer.ip}:{peer.port} chain not accepted)");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while syncing chain with {peer.ip}:{peer.port}. Error: {ex.Message}");
                }
            }

            await SyncMempoolAsync();
        }

        public async Task SyncMempoolAsync()
        {
            List<(string ip, int port)> targets;
            lock (connectedPeers)
            {
                targets = new List<(string ip, int port)>(connectedPeers);
            }

            foreach (var peer in targets)
            {
                try
                {
                    using var tcpClient = new TcpClient();
                    await tcpClient.ConnectAsync(peer.ip, peer.port);

                    using var networkStream = tcpClient.GetStream();
                    using var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    };
                    using var reader = new StreamReader(networkStream, Encoding.UTF8, leaveOpen: true);

                    var requestMessage = new NetworkMessage { Type = "GET_MEMPOOL" };
                    var jsonRequest = JsonSerializer.Serialize(requestMessage);
                    await writer.WriteLineAsync(jsonRequest);

                    var jsonResponse = await reader.ReadLineAsync();
                    if (jsonResponse == null)
                    {
                        continue;
                    }

                    var responseMessage = JsonSerializer.Deserialize<NetworkMessage>(jsonResponse);
                    if (responseMessage?.Type == "MEMPOOL")
                    {
                        var receivedTxs = responseMessage.Data.Deserialize<List<Transaction>>();
                        if (receivedTxs == null)
                        {
                            continue;
                        }

                        int addedCount = 0;
                        foreach (var tx in receivedTxs)
                        {
                            bool shouldBroadcast = false;
                            lock (chain)
                            {
                                try
                                {
                                    if (!chain.Mempool.PendingTransactions.Any(t => t.Id == tx.Id) &&
                                        !chain.Chain.SelectMany(b => b.Transactions).Any(t => t.Id == tx.Id))
                                    {
                                        chain.AddTransaction(tx);
                                        addedCount++;
                                        shouldBroadcast = true;
                                    }
                                }
                                catch (Exception ex)
                                {
                                    Console.WriteLine($"Skipped transaction {tx.Id} during mempool sync: {ex.Message}");
                                }
                            }

                            if (shouldBroadcast)
                            {
                                await BroadcastTransaction(tx);
                            }
                        }

                        Console.WriteLine($"Mempool synchronized with peer {peer.ip}:{peer.port} (added: {addedCount})");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while syncing mempool with {peer.ip}:{peer.port}. Error: {ex.Message}");
                }
            }
        }

        public async Task ListenAsync()
        {
            listener.Start();
            while (true)
            {
                try
                {
                    using var tcpClient = await listener.AcceptTcpClientAsync();
                    using var networkStream = tcpClient.GetStream();
                    using var reader = new StreamReader(networkStream, Encoding.UTF8, leaveOpen: true);

                    var jsonMessage = await reader.ReadLineAsync();
                    if (jsonMessage == null)
                    {
                        continue;
                    }

                    var message = JsonSerializer.Deserialize<NetworkMessage>(jsonMessage);
                    if (message == null)
                    {
                        continue;
                    }

                    await ProcessMessage(message, tcpClient, networkStream);
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error occurred while listening for messages. Error: {ex.Message}");
                }
            }
        }

        private async Task ProcessMessage(NetworkMessage message, TcpClient tcpClient, Stream networkStream)
        {
            switch (message.Type)
            {
                case "GET_PEERS":
                    int? requesterPort = null;
                    if (message.Data.ValueKind == JsonValueKind.Number && message.Data.TryGetInt32(out int parsedPort))
                    {
                        requesterPort = parsedPort;
                        var remoteIp = (tcpClient.Client.RemoteEndPoint as IPEndPoint)?.Address.ToString() ?? "127.0.0.1";
                        if (remoteIp == "::1" || remoteIp == IPAddress.IPv6Loopback.ToString())
                        {
                            remoteIp = "127.0.0.1";
                        }
                        AddPeer(remoteIp, parsedPort);
                    }

                    var peersList = GetKnownPeersSnapshot(requesterPort)
                        .Select(p => new PeerInfo { Ip = p.ip, Port = p.port })
                        .ToList();

                    var peersMessage = new NetworkMessage
                    {
                        Type = "PEERS",
                        Data = JsonSerializer.SerializeToElement(peersList)
                    };

                    using (var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    })
                    {
                        await writer.WriteLineAsync(JsonSerializer.Serialize(peersMessage));
                    }
                    break;

                case "TRANSACTION":
                    var tx = message.Data.Deserialize<Transaction>();
                    if (tx == null)
                    {
                        break;
                    }

                    lock (seenTransactionIds)
                    {
                        if (!seenTransactionIds.Add(tx.Id))
                        {
                            break;
                        }
                    }

                    bool addedTx = false;
                    lock (chain)
                    {
                        try
                        {
                            if (!chain.Mempool.PendingTransactions.Any(t => t.Id == tx.Id) &&
                                !chain.Chain.SelectMany(b => b.Transactions).Any(t => t.Id == tx.Id))
                            {
                                chain.AddTransaction(tx);
                                addedTx = true;
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Received invalid transaction {tx.Id}: {ex.Message}");
                        }
                    }

                    if (addedTx)
                    {
                        Console.WriteLine($"New transaction added to mempool: {tx.Id}");
                        await BroadcastTransaction(tx);
                    }
                    break;

                case "BLOCK":
                    var block = message.Data.Deserialize<Block>();
                    bool added = false;
                    if (block != null)
                    {
                        lock (chain)
                        {
                            added = chain.TryAddBlock(block);
                            if (added)
                            {
                                chain.RegisterBlockTransactionHashes(block);
                            }
                        }

                        if (!added)
                        {
                            while (true)
                            {
                                int? missingIndex = null;
                                lock (chain)
                                {
                                    var lastBlock = chain.Chain.LastOrDefault();
                                    if (lastBlock != null && block.Index > lastBlock.Index + 1)
                                    {
                                        missingIndex = lastBlock.Index + 1;
                                    }
                                }

                                if (!missingIndex.HasValue)
                                {
                                    break;
                                }

                                await RequestBlockByIndexAsync(missingIndex.Value);

                                bool recovered;
                                lock (chain)
                                {
                                    recovered = chain.GetBlockByIndex(missingIndex.Value) != null;
                                }

                                if (!recovered)
                                {
                                    break;
                                }
                            }

                            lock (chain)
                            {
                                added = chain.TryAddBlock(block);
                                if (added)
                                {
                                    chain.RegisterBlockTransactionHashes(block);
                                }
                            }
                        }
                    }

                    if (added && block != null)
                    {
                        Console.WriteLine($"New block added to the chain: {block.Index}");
                        await BroadcastBlock(block);
                    }
                    break;

                case "GET_CHAIN":
                    NetworkMessage chainMessage;
                    lock (chain)
                    {
                        chainMessage = new NetworkMessage
                        {
                            Type = "CHAIN",
                            Data = JsonSerializer.SerializeToElement(chain.Chain)
                        };
                    }

                    using (var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    })
                    {
                        await writer.WriteLineAsync(JsonSerializer.Serialize(chainMessage));
                    }
                    break;

                case "GET_MEMPOOL":
                    NetworkMessage mempoolMessage;
                    lock (chain)
                    {
                        mempoolMessage = new NetworkMessage
                        {
                            Type = "MEMPOOL",
                            Data = JsonSerializer.SerializeToElement(chain.Mempool.PendingTransactions.ToList())
                        };
                    }

                    using (var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    })
                    {
                        await writer.WriteLineAsync(JsonSerializer.Serialize(mempoolMessage));
                    }
                    break;
                case "GET_BLOCK":
                    int requestedIndex = -1;
                    if (message.Data.ValueKind == JsonValueKind.Number)
                    {
                        message.Data.TryGetInt32(out requestedIndex);
                    }

                    Block? requestedBlock;
                    lock (chain)
                    {
                        requestedBlock = chain.GetBlockByIndex(requestedIndex);
                    }

                    var blockResponse = new NetworkMessage
                    {
                        Type = requestedBlock != null ? "BLOCK" : "BLOCK_NOT_FOUND",
                        Data = JsonSerializer.SerializeToElement(requestedBlock)
                    };

                    using (var writer = new StreamWriter(networkStream, Encoding.UTF8, leaveOpen: true)
                    {
                        AutoFlush = true
                    })
                    {
                        await writer.WriteLineAsync(JsonSerializer.Serialize(blockResponse));
                    }
                    break;
                default:
                    Console.WriteLine($"Unknown message type: {message.Type}");
                    break;
            }
        }

        private class PeerInfo
        {
            public string Ip { get; set; } = string.Empty;
            public int Port { get; set; }
        }
    }
}