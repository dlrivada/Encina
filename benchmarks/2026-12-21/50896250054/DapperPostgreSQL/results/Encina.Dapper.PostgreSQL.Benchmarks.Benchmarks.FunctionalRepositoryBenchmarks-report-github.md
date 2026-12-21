```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.97 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync     | 174.3 μs | 13.75 μs | 0.75 μs |  1.06 |  15.21 KB |        1.19 |
| GetByIdAsync | 164.5 μs | 24.71 μs | 1.35 μs |  1.00 |   12.8 KB |        1.00 |
