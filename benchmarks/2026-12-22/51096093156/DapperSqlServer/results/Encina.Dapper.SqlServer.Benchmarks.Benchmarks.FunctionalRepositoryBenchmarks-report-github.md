```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 912.8 μs | 106.54 μs | 5.84 μs |  2.00 | 0.9766 |  16.58 KB |        0.90 |
| GetByIdAsync | 455.3 μs |  24.73 μs | 1.36 μs |  1.00 | 0.9766 |  18.33 KB |        1.00 |
