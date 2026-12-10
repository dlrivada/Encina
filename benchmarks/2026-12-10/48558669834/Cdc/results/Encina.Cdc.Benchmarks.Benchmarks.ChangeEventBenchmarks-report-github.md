```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.67 GB Available
.NET SDK 11.0.101
  [Host]   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method                     | Mean      | Error     | StdDev    | Ratio | Gen0   | Allocated | Alloc Ratio |
|--------------------------- |----------:|----------:|----------:|------:|-------:|----------:|------------:|
| CreateChangeEvent          | 17.880 ns | 0.4683 ns | 0.0257 ns |  0.61 | 0.0081 |     136 B |        2.43 |
| ChangeEvent_Equals         |  2.514 ns | 0.1852 ns | 0.0102 ns |  0.09 |      - |         - |        0.00 |
| ChangeEvent_WithExpression | 10.437 ns | 0.5494 ns | 0.0301 ns |  0.36 | 0.0033 |      56 B |        1.00 |
| CreateChangeMetadata       | 29.247 ns | 0.3089 ns | 0.0169 ns |  1.00 | 0.0033 |      56 B |        1.00 |
