```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.83GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.68 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 23.047 ns | 4.8962 ns | 0.2684 ns |  0.60 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  3.246 ns | 0.1839 ns | 0.0101 ns |  0.08 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 14.217 ns | 0.5705 ns | 0.0313 ns |  0.37 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 38.271 ns | 2.6973 ns | 0.1478 ns |  1.00 | 0.0033 |      56 B |        1.00 |
