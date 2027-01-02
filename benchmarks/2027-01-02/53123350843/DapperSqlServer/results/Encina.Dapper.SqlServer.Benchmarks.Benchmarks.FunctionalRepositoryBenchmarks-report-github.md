```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.24 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error        | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|-------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,583.8 μs | 10,738.95 μs | 588.64 μs |  4.56 |    1.47 |      - |  16.58 KB |        0.90 |
| GetByIdAsync |   347.2 μs |     42.61 μs |   2.34 μs |  1.00 |    0.00 | 0.9766 |  18.32 KB |        1.00 |
