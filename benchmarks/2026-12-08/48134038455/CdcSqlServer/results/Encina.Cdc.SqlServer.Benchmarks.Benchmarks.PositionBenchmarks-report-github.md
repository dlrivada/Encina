```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.25 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| ComparePositions | 2.870 ns | 0.2522 ns | 0.0138 ns |  0.50 |    0.00 |      - |         - |        0.00 |
| CreatePosition   | 5.747 ns | 0.4912 ns | 0.0269 ns |  1.00 |    0.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.302 ns | 0.7792 ns | 0.0427 ns |  1.27 |    0.01 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 7.193 ns | 3.7241 ns | 0.2041 ns |  1.25 |    0.03 | 0.0019 |      32 B |        1.33 |
