```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.17 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 342.3 μs | 1.61 μs | 2.40 μs |  1.04 | 0.4883 |  15.24 KB |        1.19 |
| GetByIdAsync | 330.5 μs | 1.91 μs | 2.85 μs |  1.00 | 0.4883 |  12.83 KB |        1.00 |
