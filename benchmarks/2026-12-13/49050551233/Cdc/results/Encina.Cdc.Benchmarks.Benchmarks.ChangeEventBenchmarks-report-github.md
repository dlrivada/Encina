```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]    : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=MediumRun  IterationCount=15  LaunchCount=2  
WarmupCount=10  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 18.504 ns | 0.0976 ns | 0.1399 ns |  0.61 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.509 ns | 0.0104 ns | 0.0149 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 11.350 ns | 0.2379 ns | 0.3335 ns |  0.38 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 30.221 ns | 0.0701 ns | 0.1005 ns |  1.00 | 0.0033 |      56 B |        1.00 |
