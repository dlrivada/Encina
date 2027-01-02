```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.5 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|----------:|------------:|
| AddAsync     | 172.5 μs | 7.95 μs | 0.44 μs |  1.12 |  15.86 KB |        1.41 |
| GetByIdAsync | 153.8 μs | 6.31 μs | 0.35 μs |  1.00 |  11.27 KB |        1.00 |
