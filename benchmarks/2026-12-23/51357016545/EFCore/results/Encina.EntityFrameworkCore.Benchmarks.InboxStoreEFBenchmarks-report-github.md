```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   355.4 μs |   425.0 μs | 23.29 μs |  1.24 |    0.22 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 8,747.4 μs | 1,249.2 μs | 68.47 μs | 30.62 |    5.11 | 2184.04 KB |       68.92 |
| AddAsync                |   156.7 μs |   362.4 μs | 19.86 μs |  0.55 |    0.11 |   23.42 KB |        0.74 |
| GetMessageAsync         |   293.3 μs | 1,089.1 μs | 59.70 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
