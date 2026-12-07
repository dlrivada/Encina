```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 9.23 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error    | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|---------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  |   840.2 μs | 336.3 μs | 18.43 μs |  1.00 |    0.00 | 0.9766 |  17.79 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 1,025.0 μs | 262.5 μs | 14.39 μs |  1.22 |    0.03 | 3.9063 |  64.07 KB |        3.60 |
