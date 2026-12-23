```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.45 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 945.7 μs | 117.28 μs | 6.43 μs |  2.06 |    0.02 | 0.9766 |  16.59 KB |        0.91 |
| GetByIdAsync | 459.6 μs |  58.68 μs | 3.22 μs |  1.00 |    0.00 | 0.9766 |  18.32 KB |        1.00 |
