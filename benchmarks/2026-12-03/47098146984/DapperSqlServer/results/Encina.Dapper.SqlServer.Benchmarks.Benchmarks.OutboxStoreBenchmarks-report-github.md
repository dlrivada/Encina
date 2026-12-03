```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.96 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean     | Error      | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |---------:|-----------:|----------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 777.7 μs | 2,900.3 μs | 158.97 μs |  1.00 |    0.00 | 0.9766 |  17.78 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 | 790.3 μs |   270.9 μs |  14.85 μs |  1.04 |    0.17 | 3.9063 |  64.04 KB |        3.60 |
