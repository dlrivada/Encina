```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.54 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error    | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|---------:|--------:|------:|----------:|------------:|
| AddAsync     | 174.7 μs | 13.63 μs | 0.75 μs |  1.11 |  15.86 KB |        1.41 |
| GetByIdAsync | 157.5 μs | 11.42 μs | 0.63 μs |  1.00 |  11.27 KB |        1.00 |
