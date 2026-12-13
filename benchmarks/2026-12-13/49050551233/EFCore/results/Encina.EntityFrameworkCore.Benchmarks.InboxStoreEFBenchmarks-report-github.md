```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.15 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  InvocationCount=1  IterationCount=15  
LaunchCount=2  UnrollFactor=1  WarmupCount=10  

```
| Method                  | Mean       | Error    | StdDev    | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|----------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   222.5 μs | 13.12 μs |  18.81 μs |  1.16 |    0.11 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,164.1 μs | 80.12 μs | 112.32 μs | 21.76 |    1.03 | 2184.04 KB |       68.92 |
| AddAsync                |   118.8 μs |  5.45 μs |   7.46 μs |  0.62 |    0.05 |   23.42 KB |        0.74 |
| GetMessageAsync         |   191.7 μs |  5.35 μs |   7.67 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
