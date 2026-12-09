```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 8.29 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean     | Error       | StdDev   | Median   | Ratio | Allocated | Alloc Ratio |
|------------------- |---------:|------------:|---------:|---------:|------:|----------:|------------:|
| BulkInsert_100Rows | 59.23 ms | 1,287.16 ms | 70.55 ms | 31.49 ms |  1.00 | 102.58 KB |        1.00 |
