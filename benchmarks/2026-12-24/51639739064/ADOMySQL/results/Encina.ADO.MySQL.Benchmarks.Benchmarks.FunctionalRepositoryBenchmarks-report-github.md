```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.84 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 750.8 μs | 132.61 μs | 7.27 μs |  2.19 |    0.02 |   6.64 KB |        1.03 |
| GetByIdAsync | 342.6 μs |  32.80 μs | 1.80 μs |  1.00 |    0.00 |   6.42 KB |        1.00 |
