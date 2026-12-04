```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 1.873 ns | 0.3061 ns | 0.0168 ns |  0.53 |    0.01 |      - |         - |        0.00 |
| CreatePosition   | 3.512 ns | 1.0056 ns | 0.0551 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 4.568 ns | 1.8595 ns | 0.1019 ns |  1.30 |    0.03 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 3.623 ns | 0.3983 ns | 0.0218 ns |  1.03 |    0.02 | 0.0019 |      32 B |        1.33 |
