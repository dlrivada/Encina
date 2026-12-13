```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 8.53 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 582.4 μs | 4.67 μs | 6.98 μs |  2.13 |    0.04 |  15.85 KB |        0.89 |
| GetByIdAsync | 273.0 μs | 2.92 μs | 4.38 μs |  1.00 |    0.00 |  17.75 KB |        1.00 |
