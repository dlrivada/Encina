```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.6 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 159.2 μs | 0.94 μs | 1.31 μs |  1.06 | 0.9766 |  15.87 KB |        1.41 |
| GetByIdAsync | 149.6 μs | 0.97 μs | 1.33 μs |  1.00 | 0.4883 |  11.29 KB |        1.00 |
