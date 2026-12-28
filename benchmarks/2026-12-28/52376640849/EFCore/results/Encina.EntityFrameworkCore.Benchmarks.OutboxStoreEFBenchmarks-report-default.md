
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.31 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

 Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
 'AddAsync single message'           |    47.45 μs |  56.50 μs |  3.097 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
 'GetPendingMessagesAsync batch=10'  |   474.44 μs | 279.08 μs | 15.297 μs | 10.03 |    0.62 |  141.82 KB |       51.14 |
 'GetPendingMessagesAsync batch=100' | 3,189.84 μs | 580.95 μs | 31.844 μs | 67.41 |    3.80 | 1297.82 KB |      467.95 |
 MarkAsProcessedAsync                |   145.10 μs | 485.15 μs | 26.592 μs |  3.07 |    0.52 |   11.71 KB |        4.22 |
