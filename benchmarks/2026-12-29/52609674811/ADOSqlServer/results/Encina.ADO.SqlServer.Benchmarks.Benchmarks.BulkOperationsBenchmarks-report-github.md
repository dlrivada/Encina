```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 7.53 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  InvocationCount=1  IterationCount=3  
LaunchCount=1  UnrollFactor=1  WarmupCount=3  

```
| Method             | Mean     | Error    | StdDev    | Ratio | Allocated | Alloc Ratio |
|------------------- |---------:|---------:|----------:|------:|----------:|------------:|
| BulkInsert_100Rows | 4.237 ms | 1.898 ms | 0.1040 ms |  1.00 |    103 KB |        1.00 |
