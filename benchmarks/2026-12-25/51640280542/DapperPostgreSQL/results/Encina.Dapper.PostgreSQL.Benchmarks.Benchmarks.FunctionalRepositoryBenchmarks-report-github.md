```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 182.4 μs | 60.65 μs | 3.32 μs |  1.09 |    0.02 | 0.7324 |  15.21 KB |        1.19 |
| GetByIdAsync | 168.1 μs | 42.61 μs | 2.34 μs |  1.00 |    0.00 | 0.7324 |   12.8 KB |        1.00 |
