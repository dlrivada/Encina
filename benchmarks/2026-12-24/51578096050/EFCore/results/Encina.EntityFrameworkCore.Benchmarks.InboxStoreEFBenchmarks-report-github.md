```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.63 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method                  | Mean       | Error      | StdDev   | Ratio | RatioSD | Allocated  | Alloc Ratio |
|------------------------ |-----------:|-----------:|---------:|------:|--------:|-----------:|------------:|
| MarkAsProcessedAsync    |   355.0 μs | 1,448.9 μs | 79.42 μs |  1.07 |    0.24 |   33.91 KB |        1.07 |
| GetExpiredMessagesAsync | 4,681.1 μs | 1,021.6 μs | 56.00 μs | 14.06 |    1.70 | 2184.04 KB |       68.92 |
| AddAsync                |   196.4 μs |   298.6 μs | 16.37 μs |  0.59 |    0.08 |   23.42 KB |        0.74 |
| GetMessageAsync         |   337.6 μs |   900.1 μs | 49.34 μs |  1.00 |    0.00 |   31.69 KB |        1.00 |
