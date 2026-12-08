```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.16 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   212.9 μs |   186.5 μs |  10.22 μs |  1.05 |    0.08 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,406.7 μs | 2,028.4 μs | 111.18 μs | 21.83 |    1.46 | 2190.35 KB |       68.85 |
| AddAsync                |   119.3 μs |   147.5 μs |   8.09 μs |  0.59 |    0.05 |   23.48 KB |        0.74 |
| GetMessageAsync         |   202.5 μs |   265.6 μs |  14.56 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
