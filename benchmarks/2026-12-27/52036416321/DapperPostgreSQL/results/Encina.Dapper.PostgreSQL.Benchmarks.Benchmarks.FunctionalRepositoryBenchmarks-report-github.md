```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.38GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 9.94 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|----------:|------------:|
| AddAsync     | 179.6 μs | 0.81 μs | 1.22 μs |  1.06 |  15.21 KB |        1.19 |
| GetByIdAsync | 168.8 μs | 0.76 μs | 1.14 μs |  1.00 |  12.81 KB |        1.00 |
