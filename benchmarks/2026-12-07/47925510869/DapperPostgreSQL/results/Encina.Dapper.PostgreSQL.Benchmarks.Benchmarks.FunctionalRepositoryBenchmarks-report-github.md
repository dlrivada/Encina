```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.77 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync     | 180.5 μs | 19.83 μs | 1.09 μs |  1.09 |  15.22 KB |        1.19 |
| GetByIdAsync | 165.9 μs |  6.91 μs | 0.38 μs |  1.00 |  12.81 KB |        1.00 |
