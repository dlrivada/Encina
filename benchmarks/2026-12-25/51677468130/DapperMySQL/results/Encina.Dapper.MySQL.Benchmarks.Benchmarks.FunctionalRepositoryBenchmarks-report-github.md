```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.63GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.7 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|--------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 751.9 μs | 7.76 μs | 11.12 μs |  2.16 |    0.04 |    8.9 KB |        1.34 |
| GetByIdAsync | 348.4 μs | 1.75 μs |  2.56 μs |  1.00 |    0.00 |   6.65 KB |        1.00 |
