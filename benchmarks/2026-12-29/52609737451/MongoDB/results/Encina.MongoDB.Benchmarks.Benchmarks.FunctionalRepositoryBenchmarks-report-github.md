```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.78GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.34 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 370.0 μs | 110.39 μs | 6.05 μs |  0.90 | 0.4883 |  20.48 KB |        0.91 |
| GetByIdAsync | 412.5 μs |  20.20 μs | 1.11 μs |  1.00 | 0.4883 |  22.42 KB |        1.00 |
