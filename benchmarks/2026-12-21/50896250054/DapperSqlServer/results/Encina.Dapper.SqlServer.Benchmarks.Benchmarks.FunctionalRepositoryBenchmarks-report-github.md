```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.39 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 855.3 μs | 2,494.55 μs | 136.73 μs |  2.52 |    0.35 | 0.9766 |  16.58 KB |        0.90 |
| GetByIdAsync | 339.5 μs |    30.38 μs |   1.67 μs |  1.00 |    0.00 | 0.9766 |  18.33 KB |        1.00 |
