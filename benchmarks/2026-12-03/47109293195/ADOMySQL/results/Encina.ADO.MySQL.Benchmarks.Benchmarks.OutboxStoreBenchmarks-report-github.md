```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.3 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                           | Mean       | Error       | StdDev   | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------------- |-----------:|------------:|---------:|------:|--------:|-------:|----------:|------------:|
| AddAsync_Single                  | 1,190.2 μs | 1,202.67 μs | 65.92 μs |  1.00 |    0.00 |      - |   6.93 KB |        1.00 |
| GetPendingMessagesAsync_Batch100 |   472.7 μs |    34.33 μs |  1.88 μs |  0.40 |    0.02 | 2.9297 |  48.64 KB |        7.02 |
