
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

 Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
 'AddAsync single message'           |    54.66 μs |  56.27 μs |  3.085 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
 'GetPendingMessagesAsync batch=10'  |   673.25 μs | 484.86 μs | 26.577 μs | 12.34 |    0.72 |  141.94 KB |       51.18 |
 'GetPendingMessagesAsync batch=100' | 4,684.72 μs | 730.09 μs | 40.019 μs | 85.89 |    4.14 | 1298.13 KB |      468.06 |
 MarkAsProcessedAsync                |   180.04 μs | 401.53 μs | 22.009 μs |  3.30 |    0.38 |   12.01 KB |        4.33 |
