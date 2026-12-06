```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.85GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.8 GB Available
.NET SDK 11.0.100
  [Host]    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method       | Mean     | Error   | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|--------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 319.6 μs | 1.54 μs | 2.25 μs |  1.04 | 0.4883 |  15.24 KB |        1.19 |
| GetByIdAsync | 306.9 μs | 1.49 μs | 2.23 μs |  1.00 | 0.4883 |  12.84 KB |        1.00 |
