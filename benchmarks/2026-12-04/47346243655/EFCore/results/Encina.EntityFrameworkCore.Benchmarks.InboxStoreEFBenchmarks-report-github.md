```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.47 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error    | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|---------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   283.6 μs | 181.7 μs |  9.96 μs |  1.15 |    0.09 |   34.03 KB |        1.07 |
| GetExpiredMessagesAsync | 8,785.6 μs | 272.0 μs | 14.91 μs | 35.52 |    2.52 | 2190.35 KB |       68.85 |
| AddAsync                |   151.9 μs | 159.4 μs |  8.74 μs |  0.61 |    0.05 |   23.48 KB |        0.74 |
| GetMessageAsync         |   248.5 μs | 371.5 μs | 20.36 μs |  1.00 |    0.00 |   31.81 KB |        1.00 |
