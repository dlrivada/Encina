
BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.26 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

 Method                              | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
------------------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
 'AddAsync single message'           |    47.14 μs |  3.206 μs |  4.599 μs |  1.00 |    0.00 |    2.77 KB |        1.00 |
 'GetPendingMessagesAsync batch=10'  |   493.16 μs | 13.247 μs | 18.570 μs | 10.55 |    1.00 |  141.82 KB |       51.14 |
 'GetPendingMessagesAsync batch=100' | 3,247.90 μs | 49.818 μs | 71.447 μs | 69.48 |    6.28 | 1298.12 KB |      468.05 |
 MarkAsProcessedAsync                |   145.00 μs |  7.546 μs | 10.328 μs |  3.10 |    0.35 |   11.71 KB |        4.22 |
