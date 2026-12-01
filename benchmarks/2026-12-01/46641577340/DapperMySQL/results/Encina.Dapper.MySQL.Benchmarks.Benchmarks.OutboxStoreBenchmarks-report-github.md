```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,927.0 μs | 31,650.06 μs | 1,734.85 μs | 1,223.3 μs |  1.00 |    0.00 |      - |    7.7 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   451.6 μs |     54.41 μs |     2.98 μs |   452.4 μs |  0.39 |    0.25 | 2.9297 |  51.19 KB |        6.65 |
