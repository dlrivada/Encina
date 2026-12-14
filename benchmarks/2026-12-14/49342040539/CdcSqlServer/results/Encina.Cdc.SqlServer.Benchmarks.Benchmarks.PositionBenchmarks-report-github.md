```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.56 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean     | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|----------------- |---------:|----------:|----------:|------:|-------:|----------:|------------:|
| ComparePositions | 2.862 ns | 0.0373 ns | 0.0020 ns |  0.46 |      - |         - |        0.00 |
| CreatePosition   | 6.180 ns | 0.2278 ns | 0.0125 ns |  1.00 | 0.0014 |      24 B |        1.00 |
| FromBytes        | 7.810 ns | 0.5248 ns | 0.0288 ns |  1.26 | 0.0014 |      24 B |        1.00 |
| ToBytes          | 6.949 ns | 1.6291 ns | 0.0893 ns |  1.12 | 0.0019 |      32 B |        1.33 |
