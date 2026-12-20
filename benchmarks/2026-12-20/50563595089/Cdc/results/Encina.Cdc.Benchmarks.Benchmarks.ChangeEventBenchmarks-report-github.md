```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| CreateChangeEvent          | 21.485 ns | 2.1698 ns | 3.2476 ns | 21.447 ns |  0.72 |    0.11 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.508 ns | 0.0098 ns | 0.0147 ns |  2.509 ns |  0.08 |    0.00 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.641 ns | 0.0980 ns | 0.1437 ns | 10.554 ns |  0.36 |    0.01 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.805 ns | 0.1708 ns | 0.2503 ns | 29.850 ns |  1.00 |    0.00 | 0.0033 |      56 B |        1.00 |
