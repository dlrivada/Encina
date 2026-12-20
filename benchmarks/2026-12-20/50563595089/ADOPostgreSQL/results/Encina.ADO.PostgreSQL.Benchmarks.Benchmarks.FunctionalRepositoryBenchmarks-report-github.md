```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.87GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.15 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|----------:|------------:|
| AddAsync     | 176.4 μs | 1.29 μs | 1.93 μs |  1.12 |  15.86 KB |        1.41 |
| GetByIdAsync | 157.4 μs | 0.63 μs | 0.94 μs |  1.00 |  11.27 KB |        1.00 |
