```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.84 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method       | Mean       | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------- |-----------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync     | 1,023.2 μs | 3,192.2 μs | 174.98 μs |  2.90 |    0.44 | 0.9766 |  16.64 KB |        0.91 |
| GetByIdAsync |   352.6 μs |   227.5 μs |  12.47 μs |  1.00 |    0.00 | 0.9766 |  18.38 KB |        1.00 |
