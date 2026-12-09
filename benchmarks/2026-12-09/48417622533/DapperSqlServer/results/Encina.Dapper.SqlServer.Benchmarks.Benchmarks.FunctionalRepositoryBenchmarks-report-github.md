```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.58 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|-------------:|------------:|-----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 3,305.9 μs | 50,259.95 μs | 2,754.92 μs | 2,096.1 μs |  9.59 |    6.92 |      - |  16.58 KB |        0.90 |
| GetByIdAsync |   344.7 μs |     24.96 μs |     1.37 μs |   344.5 μs |  1.00 |    0.00 | 0.9766 |  18.32 KB |        1.00 |
