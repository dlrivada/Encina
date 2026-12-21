```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.76GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.25 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|---------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 277.0 μs | 283.0 μs | 15.51 μs |  0.83 |    0.05 |  20.48 KB |        0.91 |
| GetByIdAsync | 336.0 μs | 205.3 μs | 11.25 μs |  1.00 |    0.00 |  22.41 KB |        1.00 |
