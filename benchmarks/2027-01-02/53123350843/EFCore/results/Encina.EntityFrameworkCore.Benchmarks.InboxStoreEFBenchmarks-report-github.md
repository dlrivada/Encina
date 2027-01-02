```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean        | Error     | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |------------:|----------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   170.25 μs | 262.21 μs | 14.373 μs |  1.05 |    0.10 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 2,196.51 μs | 594.94 μs | 32.610 μs | 13.50 |    0.81 | 2184.27 KB |       68.93 |
| AddAsync                |    98.74 μs | 180.10 μs |  9.872 μs |  0.61 |    0.06 |   23.42 KB |        0.74 |
| GetMessageAsync         |   163.20 μs | 208.41 μs | 11.423 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
