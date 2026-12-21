```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   221.1 μs | 816.7 μs | 44.77 μs |  0.84 |    0.18 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 2,543.4 μs | 430.0 μs | 23.57 μs |  9.64 |    1.17 | 2184.18 KB |       68.93 |
| AddAsync                |   124.1 μs | 444.0 μs | 24.33 μs |  0.47 |    0.10 |   23.42 KB |        0.74 |
| GetMessageAsync         |   267.2 μs | 683.5 μs | 37.46 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
