```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.05 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error     | StdDev  | Ratio | Gen0   | Allocated | Alloc Ratio |
|------------- |---------:|----------:|--------:|------:|-------:|----------:|------------:|
| AddAsync     | 313.9 μs |  22.68 μs | 1.24 μs |  0.92 | 0.9766 |  20.48 KB |        0.91 |
| GetByIdAsync | 342.1 μs | 108.79 μs | 5.96 μs |  1.00 | 0.9766 |  22.41 KB |        1.00 |
