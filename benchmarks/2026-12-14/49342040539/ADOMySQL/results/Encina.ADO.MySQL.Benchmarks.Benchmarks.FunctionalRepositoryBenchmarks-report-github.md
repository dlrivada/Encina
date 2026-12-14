```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.17 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 624.1 μs | 859.06 μs | 47.09 μs |  2.48 |    0.16 |   6.64 KB |        1.04 |
| GetByIdAsync | 251.3 μs |  53.77 μs |  2.95 μs |  1.00 |    0.00 |   6.41 KB |        1.00 |
