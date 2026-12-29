```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error       | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |-----------:|------------:|----------:|------:|--------:|----------:|------------:|
| AddAsync     | 1,019.7 μs | 6,478.83 μs | 355.13 μs |  4.09 |    1.23 |   6.64 KB |        1.03 |
| GetByIdAsync |   249.3 μs |    34.84 μs |   1.91 μs |  1.00 |    0.00 |   6.43 KB |        1.00 |
