```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.67 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|--------:|----------:|------------:|
| AddAsync     | 444.7 μs | 5.41 μs | 7.93 μs |  2.54 |    0.05 |   6.64 KB |        1.04 |
| GetByIdAsync | 175.2 μs | 0.99 μs | 1.46 μs |  1.00 |    0.00 |    6.4 KB |        1.00 |
