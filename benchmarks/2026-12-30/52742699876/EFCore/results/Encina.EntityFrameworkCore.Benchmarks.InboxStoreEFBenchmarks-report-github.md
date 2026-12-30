```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   276.2 μs |   958.9 μs | 52.56 μs |  1.23 |    0.33 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 2,649.9 μs |   736.2 μs | 40.35 μs | 11.83 |    2.51 | 2184.04 KB |       68.92 |
| AddAsync                |   152.9 μs |   272.2 μs | 14.92 μs |  0.68 |    0.16 |   23.42 KB |        0.74 |
| GetMessageAsync         |   234.1 μs | 1,127.0 μs | 61.78 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
