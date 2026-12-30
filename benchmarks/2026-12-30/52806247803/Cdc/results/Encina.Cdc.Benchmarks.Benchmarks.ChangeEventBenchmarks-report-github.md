```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 21.812 ns | 7.7356 ns | 0.4240 ns |  0.58 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.492 ns | 0.2080 ns | 0.0114 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 13.199 ns | 1.4027 ns | 0.0769 ns |  0.35 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 37.597 ns | 0.7019 ns | 0.0385 ns |  1.00 | 0.0033 |      56 B |        1.00 |
