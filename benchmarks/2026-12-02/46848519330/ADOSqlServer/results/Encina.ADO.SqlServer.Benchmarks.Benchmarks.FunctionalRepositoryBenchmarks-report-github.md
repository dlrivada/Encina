```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.99 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error        | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|-------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,782.3 μs | 15,680.60 μs | 859.51 μs |  5.20 |    2.17 | 0.9766 |  15.88 KB |        0.89 |
| GetByIdAsync |   342.6 μs |     52.41 μs |   2.87 μs |  1.00 |    0.00 | 0.9766 |  17.84 KB |        1.00 |
