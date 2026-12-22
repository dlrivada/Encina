```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.69 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error        | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|-------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,813.0 μs | 12,649.11 μs | 693.34 μs |  7.23 |    2.39 |   8.92 KB |        1.35 |
| GetByIdAsync |   250.8 μs |     40.91 μs |   2.24 μs |  1.00 |    0.00 |   6.63 KB |        1.00 |
