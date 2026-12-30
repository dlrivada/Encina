```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.38 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 420.0 μs |  39.97 μs | 2.19 μs |  0.90 | 0.9766 |  20.48 KB |        0.91 |
| GetByIdAsync | 466.0 μs | 141.03 μs | 7.73 μs |  1.00 | 0.9766 |   22.4 KB |        1.00 |
