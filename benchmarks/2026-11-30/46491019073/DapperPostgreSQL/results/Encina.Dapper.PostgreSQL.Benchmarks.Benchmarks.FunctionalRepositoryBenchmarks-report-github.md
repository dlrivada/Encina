```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.52 GB Available
.NET SDK 10.0.404
  [Host]   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  ShortRun : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync     | 187.4 μs | 22.18 μs | 1.22 μs |  1.09 |  15.16 KB |        1.19 |
| GetByIdAsync | 172.2 μs | 31.38 μs | 1.72 μs |  1.00 |  12.75 KB |        1.00 |
