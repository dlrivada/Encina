```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.64 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   314.7 μs | 805.6 μs | 44.16 μs |  1.43 |    0.23 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 4,556.2 μs | 736.9 μs | 40.39 μs | 20.74 |    2.19 | 2190.35 KB |       68.85 |
| AddAsync                |   153.1 μs | 119.7 μs |  6.56 μs |  0.70 |    0.08 |   23.48 KB |        0.74 |
| GetMessageAsync         |   222.1 μs | 530.2 μs | 29.06 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
