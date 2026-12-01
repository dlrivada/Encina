```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.52 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error     | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   218.1 μs | 124.09 μs |  6.80 μs |  1.05 |    0.12 |   34.03 KB |        1.06 |
| GetExpiredMessagesAsync | 4,210.5 μs | 406.00 μs | 22.25 μs | 20.30 |    2.18 | 2190.35 KB |       68.25 |
| AddAsync                |   118.6 μs |  52.79 μs |  2.89 μs |  0.57 |    0.06 |   23.48 KB |        0.73 |
| GetMessageAsync         |   209.4 μs | 440.97 μs | 24.17 μs |  1.00 |    0.00 |   32.09 KB |        1.00 |
