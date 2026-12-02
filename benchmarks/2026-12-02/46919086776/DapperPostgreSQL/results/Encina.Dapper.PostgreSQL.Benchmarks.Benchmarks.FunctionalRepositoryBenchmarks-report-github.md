```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.48 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync     | 177.3 μs | 20.42 μs | 1.12 μs |  1.08 |  15.22 KB |        1.19 |
| GetByIdAsync | 164.7 μs |  3.95 μs | 0.22 μs |  1.00 |  12.82 KB |        1.00 |
