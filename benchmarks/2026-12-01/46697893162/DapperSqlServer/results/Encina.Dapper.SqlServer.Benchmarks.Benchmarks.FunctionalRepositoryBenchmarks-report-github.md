```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.37GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.61 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 599.7 μs |  69.54 μs |  3.81 μs |  2.04 |    0.07 |  16.63 KB |        0.91 |
| GetByIdAsync | 294.0 μs | 214.06 μs | 11.73 μs |  1.00 |    0.00 |  18.36 KB |        1.00 |
