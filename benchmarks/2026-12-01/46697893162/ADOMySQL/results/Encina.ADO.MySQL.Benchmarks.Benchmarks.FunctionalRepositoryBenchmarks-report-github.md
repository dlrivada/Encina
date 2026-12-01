```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.34 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean     | Error        | StdDev    | Median   | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------- |---------:|-------------:|----------:|---------:|------:|--------:|----------:|------------:|
| AddAsync     | 992.7 μs | 11,872.16 μs | 650.75 μs | 622.0 μs |  3.78 |    2.15 |   6.73 KB |        1.04 |
| GetByIdAsync | 262.4 μs |     24.26 μs |   1.33 μs | 263.0 μs |  1.00 |    0.00 |   6.49 KB |        1.00 |
