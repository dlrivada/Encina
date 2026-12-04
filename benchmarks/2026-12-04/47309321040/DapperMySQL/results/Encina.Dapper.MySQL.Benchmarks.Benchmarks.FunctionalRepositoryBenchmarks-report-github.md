```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.93GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.26 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|----------:|------------:|
| AddAsync     | 734.0 μs | 108.71 μs | 5.96 μs |  2.10 |   8.96 KB |        1.34 |
| GetByIdAsync | 349.2 μs |   4.77 μs | 0.26 μs |  1.00 |   6.69 KB |        1.00 |
